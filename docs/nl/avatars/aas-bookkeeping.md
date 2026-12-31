---
title: "Synchronisatie en opslag met AAS"
description: "Welke Animator-parameters van avatars synchroniseren via Advanced Avatar Settings, het budget van 3200 bits, de verzendfrequentie, parameternamen voor menu-items, profielopslag en logregels bij synchronisatieproblemen."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "a160c41863ae"
---

Via Advanced Avatar Settings (AAS) ontvangen andere spelers de waarden van zelf toegevoegde Animator-parameters. Deze parameters synchroniseren alleen als het selectievakje Advanced Settings op [CVR Avatar](/cck/components/cvr-avatar) is aangevinkt (het vakje in de kop van het uitklapbare onderdeel Advanced Settings). Ze delen een budget van 3200 bits. Elke gesynchroniseerde float of int kost 32 bits en elke groep van maximaal acht bools kost 8 bits. Parameters die niet meer in het budget passen, blijven lokaal. Voor menu-items voor kleuren en joysticks zijn parameternamen met achtervoegsels nodig (`-r`, `-g`, `-b` en `-x`, `-y`, `-z`). Alleen parameters die bij een menu-item horen, worden in profielen opgeslagen.

## Voorwaarden voor synchronisatie [#which-parameters-sync]

Bij het laden van de avatar doorloopt het spel eenmaal de parameters van de bijbehorende `Animator` in de volgorde van de controller. Een parameter komt alleen in aanmerking voor synchronisatie als aan alle voorwaarden is voldaan. Het selectievakje Advanced Settings op CVR Avatar moet zijn aangevinkt, de naam mag niet met `#` beginnen, de parameter mag geen Trigger of [kernparameter](/avatars/animator-parameters/) zijn, mag niet door een animatiecurve worden aangestuurd en moet nog binnen het budget passen.

Het menu Advanced Settings heeft geen invloed op de selectie. Alle parameters van de controller die aan de voorwaarden voldoen, tellen mee. Ook parameters die niet meer worden gebruikt, nemen dus budget in beslag. Als Advanced Settings op een avatar is uitgeschakeld, synchroniseert geen enkele zelf toegevoegde parameter.

## Synchronisatiebudget [#bit-budget]

| Parametertype | Verbruik |
| --- | --- |
| Float | 32 bits |
| Int | 32 bits (het volledige bereik van gehele getallen wordt gesynchroniseerd) |
| Bool | 8 bits voor de eerste bool van elke groep van acht, `0` voor de volgende zeven |
| Trigger | 0 (altijd lokaal) |

Het spel controleert de parameters een voor een in de volgorde van de controller. Als het totaal door een parameter boven 3200 bits zou uitkomen, slaat het spel die over en blijft de parameter lokaal. Een latere parameter die minder bits kost, kan nog wel passen, bijvoorbeeld een bool die in een al begonnen groep valt. Houd enige ruimte in het budget, want het spel geeft geen waarschuwing als het een parameter overslaat.

De CCK toont het verbruik in het uitklapbare onderdeel Advanced Settings van CVR Avatar als `(current, generated) of 3200 Synced Bits used`. Het eerste getal geeft het verbruik van de huidige controller bij Animation Overrides aan. Het tweede geeft aan hoeveel bits de controller zou gebruiken die de CCK uit de menu-items genereert. De CCK telt ook parameters mee die door een animatiecurve worden aangestuurd. Het spel laat ze buiten beschouwing, waardoor het weergegeven verbruik iets hoger kan uitvallen dan in het spel.

## Overdracht van waarden naar andere spelers [#how-values-reach-other-players]

Andere spelers passen de waarden alleen toe als hun kopie van de avatar dezelfde gesynchroniseerde parameters heeft, met dezelfde namen en typen in dezelfde volgorde. Dat is het geval als alle clients dezelfde upload hebben geladen. Een afwijkende kopie, meestal doordat een client nog een oudere versie heeft, negeert de waarden, behoudt de standaardwaarden en schrijft de tweede logregel onder [Synchronisatieproblemen](#when-sync-fails).

De client van de speler die de avatar draagt, verzendt gewijzigde gesynchroniseerde waarden ongeveer om de vier serverticks (tien keer per seconde bij de standaardfrequentie van 40 ticks per seconde, die de server kan wijzigen). Een waarde die tussen twee verzendingen verandert en vervolgens terugkeert naar de vorige waarde, bereikt andere spelers mogelijk nooit. Een client die net waarden van die speler begint te ontvangen of een update heeft gemist, ontvangt eerst alle waarden en negeert wijzigingen totdat alle waarden binnen zijn.

Als de client van een andere speler eerder klaar is met het laden van een avatar dan de client van de speler die de avatar draagt, houdt de ontvangende client zijn kopie onzichtbaar totdat de andere client klaar is of de eerste pose en waarden zijn ontvangen. Op de componenten en scripts van de avatar worden `Awake` en `OnEnable` nog steeds uitgevoerd voordat die waarden worden toegepast. Daar zijn dus eerst de standaardwaarden uit de controller beschikbaar. Vóór 2026.4.0 activeerde de ontvanger de avatar en verborg deze vervolgens weer tijdens het wachten.

Intussen ziet die speler de [Lookalike](/avatars/lookalikes) of de vervangende figuur, met Waiting for wearer onder het naamplaatje. Een wachtende kopie vertraagt het laden van andere avatars op die client niet meer. Als de client van de speler die de avatar draagt meldt dat het laden is mislukt, bijvoorbeeld omdat een script op de avatar niet klaar is met initialiseren of omdat lokale filters de avatar blokkeren, stoppen andere spelers met het laden van hun kopie. Ze tonen dan de vervangende figuur als rood hologram met Failed to load onder het naamplaatje. Zodra de client later meldt dat de avatar is geladen, laden de andere clients de avatar opnieuw. Tijdens het downloaden meldt de client minstens elke 20 seconden de downloadvoortgang, zolang er vooruitgang is. Een trage download komt daardoor bij andere spelers niet meer over als een mislukte download.

## Parameternamen voor het menu Advanced Settings [#advanced-settings-entries-and-parameter-names]

Het spel leest elk item onder Advanced Settings uit en legt op basis van de parameternaam vast welke Animator-parameters het item aanstuurt.

| Type menu-item | Animator-parameters |
| --- | --- |
| Color | `<name>-r`, `<name>-g`, `<name>-b` |
| Joystick 3D, Input Vector 3 | `<name>-x`, `<name>-y`, `<name>-z` |
| Joystick 2D, Input Vector 2 | `<name>-x`, `<name>-y` |
| Alle overige typen (Toggle, Dropdown, Slider, Input Single) | `<name>` |

Een kleurkiezer met de naam `HairColor` heeft dus drie floatparameters op de controller nodig, namelijk `HairColor-r`, `HairColor-g` en `HairColor-b`. Een enkele parameter met de naam `HairColor` ontvangt geen waarde van de kleurkiezer. Een verwijzing vanuit een menu-item bepaalt of een parameter in een profiel kan worden opgeslagen.

## Profielopslag [#profiles]

Een profiel bewaart de waarde van elke parameter die bij een menu-item hoort, op het moment dat de speler het profiel opslaat. Kernparameters en parameters die door animatiecurven worden aangestuurd, worden niet opgeslagen. Een parameter die uitsluitend via triggers, drivers, streams of OSC wordt aangestuurd, synchroniseert wel als deze binnen het budget past, maar wordt nooit in een profiel opgeslagen.

Bij het laden van de avatar past het spel eerst de standaardwaarden van de menu-items toe en laadt vervolgens, indien aanwezig, het profiel dat de speler het laatst voor die avatar heeft geselecteerd. Bij het laden van een profiel via het menu of de OSC-aanroep `/avatar/profile/change` stelt het spel elke opgeslagen waarde op dezelfde manier in als bij het menu. De waarden synchroniseren dus net als een menuwijziging. Alleen op de lokale avatar past het spel de standaardwaarden en profielen zo toe. Andere spelers ontvangen de waarden via synchronisatie.

Het spel bewaart de profielen van elke avatar in één bestand, `<avatar id>.advavtr`, in de map `AvatarsAdvancedSettingsProfiles` binnen de gegevensmap van het spel (de map met `Player.log`, zie [Logbestanden van het spel](/logs/)). Verwijder het bestand om de standaardinstellingen van een avatar te herstellen en alle opgeslagen profielen te wissen. Een profiel onthoudt alleen de parameternamen. Na het hernoemen van een parameter stellen oude profielen die parameter niet meer in.

## Synchronisatieproblemen [#when-sync-fails]

De volgende regels in het logbestand van het spel wijzen op een probleem.

| Logregel | Betekenis |
| --- | --- |
| `Could not lay out the synced parameters of <avatar>, none of them will sync: <reason>` | De client van de speler die de avatar draagt, kon de synchronisatie-indeling niet opbouwen. Geen enkele zelf toegevoegde parameter van deze avatar synchroniseert. |
| `Ignoring <player>'s avatar settings, their copy of the avatar has different parameters from ours` | De ontvangende kopie van de avatar heeft andere gesynchroniseerde parameters, meestal omdat de twee clients verschillende versies van de avatar hebben geladen. Die kopie behoudt de standaardwaarden. |

Test de synchronisatie door op één client een menu-item te wijzigen en vanaf een tweede client in dezelfde instantie naar de avatar te kijken. Parameters die alleen op het eigen scherm veranderen, zijn lokaal. Controleer het voorvoegsel `#`, het parametertype, het budget en het selectievakje Advanced Settings op CVR Avatar. Gebruik voor deze test de geüploade avatar. Bij een Build & Test-avatar verschijnt de speler bij anderen als Incompatible (met de vervangende figuur) en verzendt het spel geen parameterwaarden (zie [Lokale builds testen](/cck/testing-and-performance#testing-local-builds)).
