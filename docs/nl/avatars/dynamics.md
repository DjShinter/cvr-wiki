---
title: "Dynamica met Dynamic Bones, Magica Cloth en wind"
description: "Secundaire beweging op avatars en props in de huidige build van het spel, met Dynamic Bones, Magica Cloth 1 en 2, onderlinge botsingen, windzones, gesynchroniseerde zwaartekracht, resets bij teleports en de contentfilters die deze systemen verwijderen."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "f9a1d757d40c"
---

Secundaire beweging omvat alles wat uit zichzelf zwaait, veert of wappert, zoals haar, staarten, oren, rokken en andere stoffen. ChilloutVR gebruikt daarvoor drie systemen, namelijk Dynamic Bones, Magica Cloth 1 en Magica Cloth 2. Deze pagina beschrijft wat het spel na het laden van een avatar of prop met deze systemen doet, van het overschrijven van cullinginstellingen en contact met de handen van andere spelers tot de invloed van wind, zwaartekracht en de contentfilters van de kijker.

## Ondersteunde systemen [#supported-systems]

Geen van de drie systemen wordt met de CCK meegeleverd. Importeer het pakket uit de Unity Asset Store in het project en gebruik de componenten zoals gebruikelijk. De CCK heeft hiervoor geen uitbreidingsmodule. Het spel heeft een eigen versie van elk systeem en voert daarmee de opgeslagen componenten uit.

| Systeem | Toegestaan op | Bijzonderheden |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | avatars, props, werelden | Het spel heeft een eigen implementatie, die op enkele punten afwijkt van de versie uit de Asset Store. Componenten met meerdere roots passen de verdelingscurven op elke root toe. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | avatars, props, werelden | Mesh cloth, bone cloth en bone spring werken alle drie. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` en de bijbehorende colliders) | avatars, props, werelden | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` en de windcomponenten van Magica Cloth 1 zijn alleen toegestaan in werelden. |
| Unity `Cloth` | alleen werelden | Het spel verwijdert deze component van avatars en props. |

Magica Cloth 2 is een apart aan te schaffen betaalde asset. Het spel verwijst ernaar met de gebruikelijke assemblynaam `MagicaClothV2`. Importeer het pakket daarom in de oorspronkelijke vorm en wijzig de naam van de assemblydefinitie niet. Raadpleeg de releaseopmerkingen voor de versie van Magica Cloth 2 die met het spel wordt meegeleverd voordat het pakket in het project wordt bijgewerkt.

## Cullinginstellingen van het spel [#culling-settings-the-game-enforces]

Bij het laden van een avatar of prop herschrijft het spel de instellingen voor cameraculling op Magica-componenten. De instellingen in de Inspector komen dus niet altijd overeen met wat in het spel wordt toegepast.

| Component | Lokale avatar | Alle andere exemplaren (avatars van andere spelers en alle props) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, mesh cloth | Cameraculling `Off` | Cameraculling `Keep` (pauzeert zolang verborgen), methode `ManualRenderer`, met de bronrenderers van de cloth als cullingrenderers |
| Magica Cloth 2, bone cloth en bone spring | Cameraculling `Off` | De ingestelde modus blijft behouden |
| Magica Cloth 1, alle cloth-typen | Het spel overschrijft de cullingmodus | Bij mesh cloth overschrijft het spel de cullingmodus, bij de overige typen blijft de ingestelde modus behouden |

De cloth-simulatie op de lokale avatar pauzeert nooit en loopt dus ook door bij het wegkijken of het gebruik van een spiegel. Als bone cloth van Magica Cloth 2 op de standaardmodus `AnimatorLinkage` staat, volgt de simulatie de `Animator` van de avatar. Het spel stelt de `Animator` van elke avatar in op Always Animate, ook bij kopieën van andere spelers. Magica vertaalt die instelling naar cullingmodus `Off`. Bone cloth op avatars van andere spelers blijft daardoor ook bewegen als geen enkele bijbehorende renderer zichtbaar is. Culling op basis van afstand, beeld en rang deactiveert nog steeds de hele avatar, inclusief cloth (zie [Schaling en culling](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)).

Op avatars schakelt het spel ook de eigen teleportafhandeling van Magica uit (in Magica Cloth 2 krijgt `teleportMode` de waarde none en in Magica Cloth 1 wordt `ResetAfterTeleport` uitgeschakeld), omdat het spel cloth zelf reset. Zie [Teleports](#teleports) hieronder.

## Botsingen tussen spelers [#intercollision]

Door onderlinge botsingen kunnen de colliders van een speler tegen Dynamic Bones en Magica Cloth 2 van andere spelers duwen. Dit gedrag hangt volledig af van de instellingen van de kijker onder Settings > Interactions > Dynamic Bone Interaction. Een avatar kan het dus niet afdwingen of uitschakelen. Magica Cloth 1 doet hier niet aan mee.

| Instelling (sleutel) | Waarden | Standaard | Functie |
|---------------|--------|---------|------------------|
| Enable Interaction (`InteractionDynamicBoneInterCollisionEnabled`) | aan, uit | aan | Hoofdschakelaar. |
| I can interact with (`InteractionDynamicBoneInterCollisionRelationFromMe`) | None, Friends, Everyone | Friends | Van wiens avatars of props de dynamica mag reageren op de colliders van de lokale speler. |
| Can interact with me (`InteractionDynamicBoneInterCollisionRelationForMe`) | None, Friends, Everyone | Friends | Wiens colliders de dynamica van de lokale speler mogen raken. |
| Global Interaction (`InteractionDynamicBoneInterCollisionRelationGlobal`) | None, Friends, Everyone | None | Botsingen tussen twee andere partijen. Bij Friends moeten beide bevriend zijn met de lokale speler. |
| Collision Placement (`InteractionDynamicBoneInterCollisionPlacement`) | Hands, HandAndFingers, Everything | Hands | Welke colliders worden gedeeld, afhankelijk van de Humanoid-bone waaronder ze staan. |

Het spel bepaalt de plaatsing van een collider door maximaal 20 niveaus omhoog te zoeken naar de dichtstbijzijnde Humanoid-bone. Hands deelt colliders onder de linker- of rechterhandbone, HandAndFingers voegt de vingerbones toe en Everything deelt alle colliders, ook die zonder bovenliggende Humanoid-bone.

Het spel beschouwt alleen de avatar van een speler als de eigen avatar of als die van een vriend. Bij props telt de vriendschapsstatus van de speler die de prop heeft gespawnd. Een zelf gespawnde prop telt daarbij noch als eigen content, noch als content van een vriend. Bij de standaardrelatie Friends raken de eigen handen dus geen cloth op zelf gespawnde props. Daarvoor is Everyone nodig.

### Standaardcolliders voor handen [#default-hand-colliders]

Om contact met de handen op elke avatar mogelijk te maken, voegt het spel bij elke Humanoid-avatar aan beide handbones een Dynamic Bone-collider en een capsulecollider van Magica Cloth 2 toe als er onder de betreffende hand nog geen collider van dat type aanwezig is. De grootte hangt af van de gemeten lengtes van de handbones. Als ergens onder een hand al een collider van dat type staat, gebruikt het spel die collider en markeert deze als handcollider. Door eigen handcolliders te plaatsen, is te bepalen hoe groot de handen zijn voor de dynamica van andere spelers.

### Gedeelde colliders [#which-colliders-are-shared]

Bij Dynamic Bones deelt het spel een collider alleen als `Bound` niet op `Inside` staat, het geen plane collider is en de grootte niet boven `0.5` uitkomt. Die grootte is de grootste aswaarde van de schaal in het wereldcoördinatenstelsel, vermenigvuldigd met de grootste waarde van de straal, de tweede straal en de hoogte. Bij Magica Cloth 2 worden plane colliders nooit gedeeld.

Plaats `NIC` tussen vierkante haken in de naam van het GameObject om een Dynamic Bone-collider alleen op de eigen content te laten werken, bijvoorbeeld `HandCollider [NIC]`. Bij de start van de collider vergelijkt het spel de naam hoofdlettergevoelig met het patroon `\[.*NIC.*\]` en schakelt bij een overeenkomst onderlinge botsingen uit voor die collider. De collider blijft dus op de eigen bones werken, maar heeft geen invloed op die van anderen. Voor colliders van Magica Cloth 2 bestaat geen dergelijk naamlabel.

### Globale botsingen voor Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Sinds 2026.4.0 gebruikt Magica Cloth 2 voor onderlinge botsingen een gedeelde pool van colliders. Voorheen werd elke toegestane collider aan elke cloth toegevoegd. Elke cloth ontvangt nu alleen colliders van avatars en props waarvan het referentiepunt binnen 3 m van het eigen referentiepunt ligt. Het spel ververst de pool ongeveer eenmaal per seconde. Zo worden haperingen in drukke instanties met Global Interaction ingeschakeld voorkomen. Voor onderlinge botsingen bij Dynamic Bones geldt geen afstandslimiet.

## Wind [#wind]

Plaats één windbron in een prop of wereld, een `WindZone` van Unity of een `MagicaWindZone` van Magica Cloth 2 (de windcomponenten van Magica Cloth 1 werken alleen in werelden). Deze werkt op alle systemen tegelijk, namelijk de eigen wind van Unity (bomen op het terrein en alles wat Unity Wind Zones uitleest), Magica Cloth 1, Magica Cloth 2 en Dynamic Bones. Bij het laden van de content voegt het spel aan dat object de bijpassende windcomponenten voor de andere systemen toe, met de instellingen uit de onderstaande tabel. Eén windbron volstaat dus. Wind uit een Magica-component zorgt er ook voor dat de wind van Unity met het object meedraait.

Windbronnen zijn alleen toegestaan op props en in werelden. Unity Wind Zones en `MagicaWindZone` zijn op avatars niet toegestaan, waardoor een avatar geen wind voor het eigen haar kan opwekken. De vroegere windinstelling voor Dynamic Bones is verdwenen. Wind heeft altijd invloed op Dynamic Bones. Met het contentfilter Wind Zones kan een kijker windzones op props verwijderen.

| Geplaatste component | Resulterende modus | Overgenomen instellingen | Niet overgenomen |
|-----------|---------|----------------------------|------------|
| Unity `WindZone`, Directional | Globale gerichte wind | Main, Turbulence, Pulse Magnitude, Pulse Frequency. De windrichting is de voorwaartse richting van het object. | |
| Unity `WindZone`, Spherical | Bolvormige radiale wind | Main, Turbulence, Pulse Magnitude, Pulse Frequency | Radius. De zone krijgt altijd een straal van `10`. Het spel stelt ook Radius op de Unity-zone zelf in op `10`. |
| `MagicaWindZone` | Dezelfde modus: global, sphere, box of sphere radial | Main, turbulentie, richtingshoeken, demping, de additieve vlag en de straal of balkafmetingen | Pulssterkte en pulsfrequentie |
| Gerichte wind van Magica Cloth 1 | Globale gerichte wind | Main, turbulentie, frequentie, richting | Pulssterkte |
| Gebiedswind van Magica Cloth 1 | Balkvormige of bolvormige gerichte wind | Main, turbulentie, frequentie, richting, straal en afmetingen van het gebied | Demping |

Voor waarden die het spel niet overneemt, gelden de standaardwaarden van het spel. De windsterkte is `5` (bereik van `0` tot `30`), turbulentie `1`, straal `10`, balkafmetingen `10` op elke as, richtingshoeken `0`, pulssterkte `0.5` en pulsfrequentie `0.5`. De dempingscurve loopt vloeiend van `1` in het midden naar `0` aan de rand en de zone is niet-additief. Dynamic Bones meten een bolvormige zone op basis van de straal maal de X-schaal van het object en een balkvormige zone in het lokale coördinatenstelsel van het object. Bij schaling van het object verandert dus ook de grootte van het gebied.

| Modus | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| Globale gerichte wind | Directional | Global | Directional wind |
| Bolvormige gerichte wind | Directional | Sphere | Area wind met de straal |
| Balkvormige gerichte wind | Directional | Box | Area wind met de balkafmetingen |
| Bolvormige radiale wind | Spherical | Sphere radial | Area wind met de straal |

### Combinatie van windzones voor Dynamic Bones [#how-dynamic-bones-combine-zones]

Dynamic Bones tellen de windkrachten op dezelfde manier op als Magica Cloth 2. Het spel meet de wind elk frame op één punt per verzameling Dynamic Bones, namelijk in het midden van de bones van de betreffende avatar of prop. Dit gebeurt dus niet per afzonderlijke bone.

1. Alle zones die op dat punt merkbare kracht uitoefenen, tellen mee. Een globale zone geldt als oneindig groot.
2. Van de niet-additieve zones levert de zone met het kleinste volume de basiskracht. Een kleine zone met windvlagen binnen een bries die door de hele wereld waait, vervangt die bries.
3. Maximaal drie additieve zones voegen hun kracht toe, in de volgorde waarin ze zijn ingeschakeld. Eventuele volgende additieve zones worden genegeerd.

## Zwaartekracht [#gravity]

Zwaartekrachtzones en wijzigingen in de zwaartekracht van de wereld beïnvloeden ook de dynamica. De richting wordt via het netwerk doorgegeven. De client van de speler neemt de op die speler toegepaste zwaartekracht op in de bewegingsgegevens. Elke andere client past die richting toe op Dynamic Bones, Magica Cloth 1 en Magica Cloth 2 van de eigen kopie van de avatar. Zo ziet iedereen het haar van de avatar in dezelfde richting vallen. Zie [Gravity Zone](/cck/components/gravity-zone) voor de zones zelf.

## Teleports [#teleports]

Bij een teleport zonder interpolatie, bijvoorbeeld bij een respawn, resetten de lokale client en alle ontvangende clients Dynamic Bones, Magica Cloth 1 en Magica Cloth 2 op de avatar met behoud van de huidige pose. Het haar en de stof springen daardoor meteen naar de nieuwe positie zonder zich over de wereld uit te rekken of te trillen. Om die reden schakelt het spel de eigen teleportdetectie van Magica op avatars uit.

## Uitschakelen van Dynamic Bones [#disabling-dynamic-bones]

Als een `DynamicBone` die het spel al simuleert wordt uitgeschakeld, bijvoorbeeld door een animatie waarmee de component of het bijbehorende GameObject wordt aan- of uitgezet, herstelt het spel de lokale positie en rotatie van de bones zoals die bij de initialisatie van de component waren. De rootbone behoudt zijn positie en krijgt alleen zijn oorspronkelijke rotatie terug als die niet in meerdere onderliggende bones vertakt. Vóór build 27541677 (2026-12-20) behielden de bones hun laatste gesimuleerde pose.

## Contentfilters [#content-filters]

De contentfilters van een kijker kunnen dynamica van een avatar of prop verwijderen voordat die verschijnt. Elk item onder Removables in Settings > Content Filters kan worden ingesteld op Hide, Friends of Show. De standaardwaarden staan in [Contentfilters](/cck/content-filtering). De tabel geeft aan wat elk filter uit de dynamicasystemen verwijdert.

| Filter | Verwijdert |
|--------|---------|
| Bone Dynamics | `DynamicBone`, bone cloth en bone spring van Magica Cloth 2 en `MagicaBoneCloth` en `MagicaBoneSpring` van Magica Cloth 1 |
| Cloth Dynamics | Mesh cloth van Magica Cloth 2, `MagicaMeshCloth` van Magica Cloth 1 |
| Bone Dynamics en Cloth Dynamics samen | `MagicaMeshSpring`, `MagicaRenderDeformer` en `MagicaVirtualDeformer` van Magica Cloth 1 |
| Dynamics Colliders | `DynamicBoneCollider`, `DynamicBonePlaneCollider` en alle colliders van Magica Cloth 1 en 2 |
| Wind Zones (alleen props) | Unity `WindZone` en `MagicaWindZone`, samen met de windcomponenten die het spel daarvoor heeft toegevoegd |

Vóór 2026.4.0 verwijderde het filter Cloth Dynamics alleen mesh cloth van Magica Cloth 2 als ook Bone Dynamics werd gefilterd. Elk filter verwijdert nu zelfstandig het bijbehorende cloth-type.

Zorg dat de avatar er ook na verwijdering van de dynamica goed uitziet. Een rok die alleen als rok herkenbaar is zolang de cloth-simulatie draait, ziet er vervormd uit voor iedereen die de dynamica wegfiltert. Stel ter controle Bone Dynamics en Cloth Dynamics in op Hide en laat Filter Own Avatar ingeschakeld (deze instelling past de filters toe op de eigen avatar en staat standaard aan). Herlaad de avatar en bekijk deze in een spiegel.

## Verwante onderwerpen [#related]

[Schaling en culling](/avatars/scaling-and-culling) beschrijft wat er met dynamica gebeurt als culling avatars van andere spelers verbergt. [CVR Avatar](/cck/components/cvr-avatar) is de hoofdcomponent en [CVR Pointer](/cck/components/cvr-pointer) legt uit waarom pointers niet onder Magica Cloth horen.
