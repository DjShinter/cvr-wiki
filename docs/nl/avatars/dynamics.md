---
title: "Dynamica met Dynamic Bones, Magica Cloth en wind"
description: "Secundaire beweging op avatars en props, met Dynamic Bones, Magica Cloth 1 en 2, onderlinge botsingen, het CVRWindZone-windsysteem, gesynchroniseerde zwaartekracht, teleports en contentfilters."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "40a9c2c6f8bf"
---

Secundaire beweging is de vrije beweging van bijvoorbeeld haar, staarten, oren, rokken en andere stoffen. ChilloutVR ondersteunt hiervoor Dynamic Bones, Magica Cloth 1 en Magica Cloth 2 en bepaalt bij het laden van een avatar of prop hoe culling, contact met andere spelers, wind, zwaartekracht en contentfilters op deze systemen worden toegepast.

## Ondersteunde systemen [#supported-systems]

Deze drie systemen worden los van de CCK geleverd en hebben geen extra CCK-module nodig. Importeer het pakket uit de Unity Asset Store en gebruik de componenten zoals gebruikelijk. Het spel voert de geserialiseerde componenten uit met de eigen versie van elk systeem.

| Systeem | Toegestaan op | Bijzonderheden |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | avatars, props, werelden | Het spel gebruikt een eigen implementatie op basis van jobs (`Zettai.DbJobsAvatarManager`). Componenten met meerdere roots passen hun verdelingscurven toe op elke root. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | avatars, props, werelden | Werkt zonder CCK-module. Mesh cloth, bone cloth en bone spring worden alle ondersteund. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` en de bijbehorende colliders) | avatars, props, werelden | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` en de windcomponenten van Magica Cloth 1 zijn alleen toegestaan in werelden. |
| Unity `Cloth` | alleen werelden | Het spel verwijdert deze component van avatars en props. |

Magica Cloth 2 is een apart verkrijgbaar betaald pakket. Het spel verwijst ernaar via de gebruikelijke assemblynaam `MagicaClothV2`. Importeer het pakket daarom zonder de assemblydefinitie te hernoemen. De huidige spelbuild legt niet vast welke versie van Magica Cloth 2 is meegeleverd. Raadpleeg de releaseopmerkingen voordat het pakket in een project wordt bijgewerkt.

## Cullinginstellingen van het spel [#culling-settings-the-game-enforces]

Wanneer een avatar of prop laadt, kan het spel de instellingen voor cameraculling van Magica-componenten uit de Inspector overschrijven.

| Component | Lokale avatar | Alle andere exemplaren (avatars van andere spelers en alle props) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, mesh cloth | Cameraculling `Off` | Cameraculling `Keep` (pauzeert zolang verborgen), methode `ManualRenderer` met de eigen bronrenderers als cullingrenderers |
| Magica Cloth 2, bone cloth en bone spring | Cameraculling `Off` | De ingestelde modus blijft behouden |
| Magica Cloth 1, alle cloth | Cullingmodus wordt overschreven | Bij mesh cloth wordt de modus overschreven, bij de overige typen blijft de ingestelde modus behouden |

Op de lokale avatar blijft de cloth-simulatie altijd draaien, ook bij wegkijken of in een spiegel. In de standaardmodus `AnimatorLinkage` volgt bone cloth van Magica Cloth 2 de `Animator` van de avatar. Bij andere spelers stelt het spel de Animator in op Cull Update Transforms. Dat correspondeert met `Reset`, waardoor bone cloth op die avatars wordt gereset zodra geen van de bijbehorende renderers zichtbaar is.

Voor avatars schakelt het spel de teleportafhandeling van Magica zelf uit. In Magica Cloth 2 krijgt `teleportMode` de waarde none en in Magica Cloth 1 schakelt het spel `ResetAfterTeleport` uit. Het spel verzorgt de reset zelf, zoals beschreven onder [Teleports](#teleports).

## Botsingen tussen spelers [#intercollision]

Met onderlinge botsingen kunnen de colliders van een speler invloed uitoefenen op Dynamic Bones en Magica Cloth 2 van een andere speler. `CVRDynamicsManager` voert dit uit volgens de instellingen van de kijker. Een avatar kan dit gedrag niet afdwingen of uitschakelen. Magica Cloth 1 doet niet mee.

| Instellingssleutel | Waarden | Waarde na migratie van instellingen | Functie |
|-------------|--------|-------------------------------------|------------------|
| `InteractionDynamicBoneInterCollisionEnabled` | aan, uit | aan | Hoofdschakelaar. |
| `InteractionDynamicBoneInterCollisionRelationFromMe` | `None`, `Friends`, `Everyone` | `Friends` | Van wie de dynamica op colliders van de lokale speler mag reageren. |
| `InteractionDynamicBoneInterCollisionRelationForMe` | `None`, `Friends`, `Everyone` | `Friends` | Wiens colliders de dynamica van de lokale speler mogen raken. |
| `InteractionDynamicBoneInterCollisionRelationGlobal` | `None`, `Friends`, `Everyone` | `None` | Botsingen tussen twee andere partijen. Bij `Friends` moeten beide bevriend zijn met de lokale speler. |
| `InteractionDynamicBoneInterCollisionPlacement` | `Hands`, `HandAndFingers`, `Everything` | `Hands` | Welke colliders worden gedeeld, op basis van de bovenliggende Humanoid-bone. |

Voor de plaatsing van een collider zoekt het spel maximaal 20 niveaus omhoog naar de dichtstbijzijnde Humanoid-bone. `Hands` deelt colliders onder de linker- of rechterhandbone en `HandAndFingers` voegt de vingerbones toe. `Everything` deelt alle colliders, ook zonder bovenliggende Humanoid-bone.

Het spel behandelt alleen de avatar van een speler als de eigen avatar of als die van een vriend. Voor props telt de vriendschapsstatus van de speler die de prop heeft gespawnd. Een zelf gespawnde prop valt buiten beide categorieën. Met de standaardrelatie `Friends` raken de eigen handen daardoor geen cloth op zelf gespawnde props. Daarvoor is `Everyone` nodig.

### Standaardcolliders voor handen [#default-hand-colliders]

Op elke handbone van een Humanoid-avatar voegt het spel een Dynamic Bone-collider en een Magica Cloth 2-capsulecollider toe als er onder die hand nog geen collider van het betreffende type staat. De lengte van de handbones bepaalt de grootte. Als er al een collider van dat type onder de hand staat, gebruikt en markeert het spel die als handcollider. Plaats eigen handcolliders om te bepalen hoe groot de handen zijn voor de dynamica van andere spelers.

### Gedeelde colliders [#which-colliders-are-shared]

Bij Dynamic Bones slaat het spel een collider over als `Bound` op `Inside` staat, als het een plane collider is of als de grootte meer dan `0.5` bedraagt. De grootte is de grootste aswaarde van de wereldschaal maal de grootste waarde van straal, tweede straal en hoogte. Bij Magica Cloth 2 worden plane colliders nooit gedeeld.

Plaats `NIC` tussen vierkante haken in de naam van het GameObject om een Dynamic Bone-collider lokaal te houden, bijvoorbeeld `HandCollider [NIC]`. Bij de start van de collider vergelijkt het spel de naam hoofdlettergevoelig met `\[.*NIC.*\]`. Bij een overeenkomst schakelt het onderlinge botsingen voor die collider uit. De collider blijft op de eigen bones werken. Voor colliders van Magica Cloth 2 bestaat geen overeenkomstige naamtag.

### Globale botsingen voor Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Vanaf 2026.4.0 gebruikt Magica Cloth 2 voor onderlinge botsingen een gedeelde pool van colliders. Elke cloth ontvangt alleen colliders van avatars en props waarvan het referentiepunt binnen 3 m van het eigen referentiepunt ligt. Het spel ververst de pool ongeveer eenmaal per seconde. Dit voorkomt haperingen in drukke instanties met globale botsingen ingeschakeld. Voor Dynamic Bones geldt deze afstandsgrens niet.

## Wind [#wind]

Alle wind in het spel loopt via `ABI.CCK.Components.CVRWindZone` in `Assembly-CSharp.dll`. Deze component ontbreekt in de CCK. Tijdens het laden van een wereld of prop plaatst het spel een `CVRWindZone` naast elke Unity-`WindZone`, Magica Cloth 2-`MagicaWindZone` en windcomponent van Magica Cloth 1. Het neemt de instellingen over en maakt de ontbrekende equivalenten op hetzelfde object aan. Eén zone stuurt zo Unity-wind (voor terreinbomen en andere onderdelen die Unity Wind Zones uitlezen), Magica Cloth 1, Magica Cloth 2 en Dynamic Bones tegelijk aan.

Windbronnen zijn uitsluitend toegestaan op props en in werelden. Op avatars zijn Unity Wind Zones, `MagicaWindZone` en `CVRWindZone` niet toegestaan. Een avatar kan dus geen wind voor het eigen haar opwekken. De oude windinstelling voor Dynamic Bones is verdwenen. Wind werkt altijd op Dynamic Bones. Met het contentfilter voor windzones kan de kijker windzones op props verwijderen.

| Veld van `CVRWindZone` | Standaard | Bereik | Bijzonderheden |
|---------------------|---------|-------|-------|
| `mode` | `GlobalDirectional` | | Zie de modi hieronder. |
| `windMain` | `5` | `0` tot `30` | Sterkte. |
| `windTurbulence` | `1` | `0` tot `1` | |
| `radius` | `10` | | Bolvormige modi. |
| `boxSize` | `(10, 10, 10)` | | Balkvormige modus. |
| `directionAngleX`, `directionAngleY` | `0` | `-180` tot `180` | Richting voor de gerichte modi, relatief aan het object. |
| `windPulseMagnitude` | `0.5` | `0` tot `1` | Wordt doorgegeven aan de wind van Unity. |
| `windPulseFrequency` | `0.5` | `0` tot `10` | Wordt doorgegeven aan de wind van Unity en Magica Cloth 1. |
| `attenuation` | vloeiend van `1` naar `0` | | Afname van het midden naar de rand van het gebied. |
| `isAddition` | `false` | | Additieve zone, zoals hieronder beschreven. |

| Modus | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| `GlobalDirectional` | Directional | Global | `MagicaDirectionalWind` |
| `SphereDirectional` | Directional | Sphere | `MagicaAreaWind` met `radius` |
| `BoxDirectional` | Directional | Box | `MagicaAreaWind` met `boxSize` |
| `SphereRadial` | Spherical | Sphere radial | `MagicaAreaWind` met `radius` |

Bij omzetting wordt een Unity Wind Zone in de modus Directional een `GlobalDirectional` en een zone in Spherical een `SphereRadial`, met behoud van sterkte, turbulentie en beide pulswaarden. Een `MagicaWindZone` behoudt de modus, sterkte, turbulentie, richting, afnamecurve, grootte en additieve vlag. Een gerichte windcomponent in Magica Cloth 1 wordt `GlobalDirectional` en een gebiedscomponent `BoxDirectional` of `SphereDirectional`. Velden die in de bron ontbreken, behouden de standaardwaarden hierboven.

### Combinatie van windzones voor Dynamic Bones [#how-dynamic-bones-combine-zones]

Dynamic Bones combineren wind op dezelfde manier als Magica Cloth 2. Het spel meet de wind elk frame op één punt per verzameling Dynamic Bones, in het midden van de bones van de avatar of prop.

1. Alle zones die op dat punt merkbare kracht uitoefenen, tellen mee. Een globale zone geldt als oneindig groot.
2. Van de niet-additieve zones levert die met het kleinste volume de basiskracht. Een kleine zone met windvlagen binnen een wereldwijde bries vervangt dus die bries.
3. Maximaal drie additieve zones voegen hun kracht toe, in de volgorde waarin ze zijn ingeschakeld. Overige additieve zones tellen niet mee.

## Zwaartekracht [#gravity]

Zwaartekrachtzones en gewijzigde wereldzwaartekracht beïnvloeden ook de dynamica. De lokale client neemt de toegepaste zwaartekrachtrichting op in het bewegingspakket. Andere clients passen die richting toe op Dynamic Bones, Magica Cloth 1 en Magica Cloth 2 op hun kopie van de avatar. De clients hoeven zwaartekracht dus niet afzonderlijk voor elke avatar in de instantie te bepalen en tonen het haar voor iedereen in dezelfde richting. Zie [Gravity Zone](/cck/components/gravity-zone) voor de zones zelf.

## Teleports [#teleports]

Bij een teleport zonder interpolatie, bijvoorbeeld bij een respawn, verhoogt de lokale client een continuïteitsteller die meegaat in het bewegingspakket. De lokale client en alle ontvangende clients resetten dan Dynamic Bones, Magica Cloth 1 en Magica Cloth 2 op de avatar met behoud van de huidige pose. Haar en stof springen daardoor meteen naar de nieuwe positie zonder uit te rekken of te trillen. Daarom schakelt het spel Magica’s eigen teleportdetectie op avatars uit.

## Contentfilters [#content-filters]

De contentfilters van de kijker kunnen dynamica van een avatar of prop verwijderen voordat die verschijnt. De pagina [Contentfilters](/cck/content-filtering) beschrijft de filters en standaardwaarden. De onderstaande tabel toont wat elk filter uit de dynamicasystemen verwijdert.

| `Removable`-vlag | Verwijdert |
|------------------|---------|
| `DynamicBones` | `DynamicBone`, bone cloth en bone spring van Magica Cloth 2, en `MagicaBoneCloth` en `MagicaBoneSpring` van Magica Cloth 1 |
| `DynamicMesh` | Mesh cloth van Magica Cloth 2 en `MagicaMeshCloth` van Magica Cloth 1 |
| `DynamicBones` en `DynamicMesh` samen | `MagicaMeshSpring`, `MagicaRenderDeformer` en `MagicaVirtualDeformer` van Magica Cloth 1 |
| `DynamicsColliders` | `DynamicBoneCollider`, `DynamicBonePlaneCollider` en alle colliders van Magica Cloth 1 en 2 |
| `WindZone` | Unity-`WindZone`, `MagicaWindZone` en `CVRWindZone` op props |

Vóór 2026.4.0 verwijderde het filter Dynamic Mesh alleen mesh cloth van Magica Cloth 2 als ook Dynamic Bones werd gefilterd. Elk filter verwijdert nu zelfstandig het bijbehorende cloth-type.

Zorg dat de avatar er ook zonder dynamica goed uitziet. Een rok die alleen door de cloth-simulatie zijn vorm krijgt, ziet er verkeerd uit voor kijkers die deze simulatie wegfilteren.

## Verwante onderwerpen [#related]

[Schaling en culling](/avatars/scaling-and-culling) beschrijft wat er met dynamica gebeurt bij culling van avatars van andere spelers. [CVR Avatar](/cck/components/cvr-avatar) is de hoofdcomponent van de avatar. [CVR Pointer](/cck/components/cvr-pointer) beschrijft waarom pointers niet onder Magica Cloth horen.
