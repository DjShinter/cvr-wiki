---
title: "Dynamik med Dynamic Bones, Magica Cloth og vind"
description: "Det aktuelle klientbuilds simulering af sekundær bevægelse på avatarer og props med Dynamic Bones, Magica Cloth 1 og 2, kollisioner mellem spilleres dynamikkomponenter, vindzoner, netværkssynkroniseret tyngdekraft, nulstilling ved teleportering og indholdsfiltre."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "f9a1d757d40c"
---

Sekundær bevægelse er de bevægelser, der opstår, når f.eks. hår, haler, ører, skørter og andet stof svajer, hopper eller bølger af sig selv. ChilloutVR bruger tre systemer til at simulere dem: Dynamic Bones, Magica Cloth 1 og Magica Cloth 2. Efter indlæsning af en avatar eller prop styrer spillet, hvilke indstillinger for frasortering der overskrives, hvordan andre spilleres hænder påvirker dynamikkomponenterne, hvordan vind og tyngdekraft virker på dem, og hvad andre spilleres indholdsfiltre fjerner.

## Understøttede systemer [#supported-systems]

Ingen af de tre systemer følger med CCK. Importér pakken fra Unity Asset Store i dit projekt, og brug komponenterne som normalt. CCK har intet tilføjelsesmodul til dem. Spillet bruger sin egen kopi af hvert system til at køre de gemte komponenter.

| System | Tilladt indhold | Bemærkninger |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | avatarer, props, verdener | Spillet bruger sin egen implementering, så enkelte detaljer afviger fra versionen i Asset Store. Komponenter med flere rødder anvender fordelingskurverne på hver rod. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | avatarer, props, verdener | Mesh cloth, bone cloth og bone spring fungerer alle. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` og tilhørende collidere) | avatarer, props, verdener | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` og vindkomponenterne fra Magica Cloth 1 er kun tilladt i verdener. |
| Unity `Cloth` | kun verdener | Spillet fjerner komponenten fra avatarer og props. |

Magica Cloth 2 er et asset, der købes separat. Spillet henviser til det via det sædvanlige assemblynavn `MagicaClothV2`, så importér pakken som leveret, og behold navnet på dens assemblydefinition. Kontrollér i udgivelsesnoterne, hvilken version af Magica Cloth 2 der følger med spillet, inden du opgraderer pakken i projektet.

## Spillets indstillinger for frasortering [#culling-settings-the-game-enforces]

Når en avatar eller prop indlæses, overskriver spillet indstillingerne for kamerabaseret frasortering på Magica-komponenter. Indstillingerne i Inspector gælder derfor ikke altid i spillet.

| Komponent | Din egen avatar | Alle andre kopier (andre spilleres avatarer og alle props) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, mesh cloth | Kamerabaseret frasortering på `Off` | Kamerabaseret frasortering på `Keep` (pause, mens objektet er skjult), metoden `ManualRenderer` og stoffets egne kilderenderere som grundlag for frasorteringen |
| Magica Cloth 2, bone cloth og bone spring | Kamerabaseret frasortering på `Off` | Spillet bevarer din indstilling |
| Magica Cloth 1, alle stoftyper | Spillet overskriver frasorteringstilstanden | Spillet overskriver frasorteringstilstanden for mesh cloth og bevarer din indstilling for øvrige stoftyper |

Stofsimuleringen på din egen avatar sættes aldrig på pause, så den fortsætter, mens du kigger væk eller bruger et spejl. Hvis du beholder standardtilstanden `AnimatorLinkage` for bone cloth i Magica Cloth 2, følger frasorteringen avatarens `Animator`. Spillet sætter alle avatarers `Animator` til Always Animate, også på kopier af andre spilleres avatarer. Magica omsætter denne indstilling til frasorteringstilstanden `Off`, så bone cloth på andre spilleres avatarer stadig simuleres, selv om ingen af dens renderere er synlige. Frasortering efter afstand, synsfelt og rang deaktiverer dog stadig hele avataren, inklusive stoffet (se [Skalering og frasortering](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)).

På avatarer slår spillet også Magicas egen håndtering af teleportering fra. I Magica Cloth 2 sættes `teleportMode` til none, og i Magica Cloth 1 slås `ResetAfterTeleport` fra, fordi spillet selv nulstiller stoffet. Se [Teleportering](#teleports) nedenfor.

## Kollision mellem spilleres dynamikkomponenter [#intercollision]

Med denne funktion kan én spillers collidere skubbe til en anden spillers Dynamic Bones og Magica Cloth 2. Funktionen styres udelukkende af indstillingerne hos hver spiller, der ser avataren, under Settings > Interactions > Dynamic Bone Interaction. Du kan derfor ikke tvinge funktionen til eller fra via din avatar. Magica Cloth 1 deltager ikke.

| Indstilling (nøgle) | Værdier | Standard | Virkning |
|---------------|--------|---------|------------------|
| Enable Interaction (`InteractionDynamicBoneInterCollisionEnabled`) | til, fra | til | Slår hele funktionen til eller fra. |
| I can interact with (`InteractionDynamicBoneInterCollisionRelationFromMe`) | None, Friends, Everyone | Friends | Hvilke spilleres dynamikkomponenter dine collidere må påvirke. |
| Can interact with me (`InteractionDynamicBoneInterCollisionRelationForMe`) | None, Friends, Everyone | Friends | Hvilke spilleres collidere der må påvirke dine dynamikkomponenter. |
| Global Interaction (`InteractionDynamicBoneInterCollisionRelationGlobal`) | None, Friends, Everyone | None | Kollisioner mellem to andre parter. Med Friends skal begge være dine venner. |
| Collision Placement (`InteractionDynamicBoneInterCollisionPlacement`) | Hands, HandAndFingers, Everything | Hands | Hvilke collidere der deles, ud fra den knogle i Humanoid-rigget, de sidder under. |

Spillet bestemmer colliderens placering ved at søge op gennem dens overordnede objekter efter den nærmeste Humanoid-knogle (højst 20 niveauer). Hands deler collidere under venstre eller højre håndknogle, HandAndFingers medtager fingerknoglerne, og Everything deler samtlige collidere, også dem, der ikke sidder under nogen Humanoid-knogle.

Kun spilleravatarer kan tælle som din egen avatar eller som en vens avatar. For props gælder vennestatus for den spiller, der spawnede proppen. En prop, du selv har spawnet, tæller hverken som din egen avatar eller som en vens. Med standardindstillingen Friends påvirker dine hænder derfor ikke stoffet på dine egne props. Det kræver Everyone.

### Standardcollidere til hænder [#default-hand-colliders]

For at hænderne fungerer på alle Humanoid-avatarer, tilføjer spillet en Dynamic Bone-collider og en Magica Cloth 2-kapselcollider på hver håndknogle, hvis der ikke allerede findes en collider af den pågældende type under hånden. Størrelsen beregnes ud fra håndens målte knoglelængder. Hvis der allerede findes en collider af den pågældende type et sted under hånden, markerer spillet den som håndcollider og bruger den. Ved at placere dine egne håndcollidere kan du styre størrelsen af det område, hvor hænderne påvirker andre spilleres dynamikkomponenter.

### Delte collidere [#which-colliders-are-shared]

Kun visse collidere deltager i kollisioner mellem spillere. For Dynamic Bones springes en collider over, hvis dens `Bound` er `Inside`, hvis den er plan, eller hvis dens størrelse overstiger `0.5`. Størrelsen er produktet af den største komponent i objektets skalering i verdenskoordinater og den største af radius, sekundær radius og højde. Magica Cloth 2 deler aldrig plane collidere.

Sæt `NIC` i kantede parenteser i navnet på colliderens GameObject, f.eks. `HandCollider [NIC]`, hvis en Dynamic Bone-collider skal holdes lokal. Når collideren starter, søger spillet efter mønsteret `\[.*NIC.*\]` med forskel på store og små bogstaver. Finder det mønsteret, slår det kollision mellem spilleres dynamikkomponenter fra for collideren, så den stadig påvirker dine egne knogler, men ingen andres. Magica Cloth 2-collidere har ingen tilsvarende navnemarkør.

### Globale kollisioner i Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Siden 2026.4.0 bruger Magica Cloth 2 en fælles pulje af collidere til kollisioner mellem spilleres dynamikkomponenter, så hver stofkomponent ikke længere får tilføjet alle tilladte collidere. En stofkomponent modtager kun collidere fra avatarer og props, hvis referencepunkt ligger inden for 3 m af dens eget referencepunkt. Spillet opdaterer puljen omtrent én gang i sekundet. Det forhindrer hak i spillet i fyldte instanser med Global Interaction slået til. Kollisioner mellem spilleres Dynamic Bones har ingen tilsvarende afstandsgrænse.

## Vind [#wind]

Placér én vindkilde på en prop eller i en verden, enten en Unity `WindZone` eller en `MagicaWindZone` fra Magica Cloth 2 (vindkomponenterne fra Magica Cloth 1 fungerer kun i verdener). Vinden påvirker alle systemerne: Unitys egen vind til terrænets træer og alt andet, der bruger Unity Wind Zones, samt Magica Cloth 1, Magica Cloth 2 og Dynamic Bones. Når indholdet indlæses, tilføjer spillet de tilsvarende vindkilder til de øvrige systemer på samme objekt med indstillingerne i tabellen nedenfor. Én vindkilde er derfor tilstrækkelig. En vindkilde fra Magica får også Unitys vindretning til at følge objektets rotation.

Vindkilder er kun tilladt på props og i verdener. Unity Wind Zone og `MagicaWindZone` er ikke tilladt på avatarer, så en avatar kan ikke skabe vind i sit eget hår. Den tidligere vindindstilling for Dynamic Bones er fjernet. Vind påvirker altid Dynamic Bones, og spillere, der ikke ønsker det, kan fjerne vindzoner fra props med indholdsfilteret Wind Zones.

| Placeret komponent | Resulterende tilstand | Kopierede indstillinger | Indstillinger, der ikke kopieres |
|-----------|---------|----------------------------|------------|
| Unity `WindZone`, Directional | Global vind med fast retning | Main, Turbulence, Pulse Magnitude, Pulse Frequency. Retningen svarer til objektets fremadvektor. | |
| Unity `WindZone`, Spherical | Radial vind i en kugle | Main, Turbulence, Pulse Magnitude, Pulse Frequency | Radius. Zonen får altid radius `10`, og spillet sætter også Radius på Unitys egen zone til `10`. |
| `MagicaWindZone` | Samme tilstand: global, sphere, box eller sphere radial | Main, turbulens, retningsvinkler, dæmpning, indstillingen for additiv vind og radius eller kassestørrelse | Pulsens styrke og frekvens |
| Retningsbestemt vind fra Magica Cloth 1 | Global vind med fast retning | Main, turbulens, frekvens, retning | Pulsens styrke |
| Områdevind fra Magica Cloth 1 | Vind med fast retning i en kasse eller kugle | Main, turbulens, frekvens, retning, områdets radius og størrelse | Dæmpning |

Værdier, der ikke kopieres, beholder spillets standardværdier: styrke `5` (interval fra `0` til `30`), turbulens `1`, radius `10`, kassestørrelse `10` på hver akse, retningsvinkler `0`, pulsstyrke `0.5`, pulsfrekvens `0.5`, en dæmpningskurve med blød overgang fra `1` i centrum til `0` ved kanten og ingen additiv vind. Dynamic Bones beregner en kuglezones størrelse som radius ganget med objektets skalering langs X-aksen og måler en kassezone i objektets lokale koordinater. Når objektet skaleres, skaleres området derfor også.

| Tilstand | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| Global vind med fast retning | Directional | Global | Retningsbestemt vind |
| Vind med fast retning i en kugle | Directional | Sphere | Områdevind med den angivne radius |
| Vind med fast retning i en kasse | Directional | Box | Områdevind med den angivne kassestørrelse |
| Radial vind i en kugle | Spherical | Sphere radial | Områdevind med den angivne radius |

### Kombination af vindzoner i Dynamic Bones [#how-dynamic-bones-combine-zones]

Dynamic Bones kombinerer vind på samme måde som Magica Cloth 2. For hvert billede måler spillet vinden ét sted pr. sæt Dynamic Bones (i centrum af avatarens eller proppens knogler). Vinden måles altså ikke særskilt for hver knogle.

1. Spillet medtager alle zoner, der giver en mærkbar kraft i punktet. En global zone regnes som uendeligt stor.
2. Af zonerne uden additiv vind leverer den med det mindste volumen grundkraften. En lille zone med vindstød i en verden med en gennemgående brise erstatter derfor brisen.
3. Spillet lægger kraften fra op til tre additive zoner til i den rækkefølge, de blev aktiveret. Øvrige additive zoner ignoreres.

## Tyngdekraft [#gravity]

Tyngdekraftszoner og ændringer i verdens tyngdekraft påvirker også dynamikkomponenternes bevægelse. Retningen synkroniseres over netværket. Din klient føjer retningen af den tyngdekraft, der påvirker dig, til dine bevægelsesdata. Alle andre klienter anvender retningen på Dynamic Bones, Magica Cloth 1 og Magica Cloth 2 på deres kopi af din avatar, så alle ser dit hår falde i samme retning. Se [Gravity Zone](/cck/components/gravity-zone) for selve zonerne.

## Teleportering [#teleports]

Når du teleporterer uden interpolation, f.eks. ved respawn, nulstiller både din egen og alle andre klienter Dynamic Bones, Magica Cloth 1 og Magica Cloth 2 på din avatar, mens deres aktuelle positur bevares. Hår og stof følger dermed direkte med til den nye position uden at strække sig hen over verdenen eller ryste. Derfor slår spillet Magicas egen registrering af teleportering fra på avatarer.

## Deaktivering af Dynamic Bones [#disabling-dynamic-bones]

Når en `DynamicBone`, som spillet allerede simulerer, deaktiveres, f.eks. af en animation, der slår komponenten eller dens GameObject fra, fører spillet knoglerne tilbage til den lokale position og rotation, de havde ved komponentens opsætning. Rodknoglen beholder sin position og får kun sin oprindelige rotation tilbage, hvis den ikke forgrener sig i flere underordnede knogler. Før build 27541677 (2026-12-20) beholdt knoglerne deres senest simulerede positur.

## Indholdsfiltre [#content-filters]

En anden spillers indholdsfilter kan fjerne dynamikkomponenter fra din avatar eller prop, inden den vises. Hver indstilling under Removables i Settings > Content Filters kan sættes til Hide, Friends eller Show. [Indholdsfiltrering](/cck/content-filtering) angiver standardværdierne. Tabellen viser, hvilke dele af dynamiksystemerne hvert filter fjerner.

| Filter | Fjerner |
|--------|---------|
| Bone Dynamics | `DynamicBone`, bone cloth og bone spring fra Magica Cloth 2 samt `MagicaBoneCloth` og `MagicaBoneSpring` fra Magica Cloth 1 |
| Cloth Dynamics | Mesh cloth fra Magica Cloth 2 og `MagicaMeshCloth` fra Magica Cloth 1 |
| Bone Dynamics og Cloth Dynamics sammen | `MagicaMeshSpring`, `MagicaRenderDeformer` og `MagicaVirtualDeformer` fra Magica Cloth 1 |
| Dynamics Colliders | `DynamicBoneCollider`, `DynamicBonePlaneCollider` og alle collidere fra Magica Cloth 1 og 2 |
| Wind Zones (kun props) | Unity `WindZone` og `MagicaWindZone` samt de tilsvarende vindkilder, spillet har tilføjet |

Før 2026.4.0 fjernede filteret Cloth Dynamics kun mesh cloth fra Magica Cloth 2, hvis Bone Dynamics også var filtreret fra. Nu fjerner hvert filter sin egen stoftype uafhængigt af det andet.

Byg din avatar, så den stadig ser rigtig ud efter fjernelse af dynamikkomponenterne. Et skørt, der kun ligner et skørt under stofsimulering, ser forkert ud for alle, der filtrerer den fra. Sæt Bone Dynamics og Cloth Dynamics til Hide for at kontrollere dette. Lad Filter Own Avatar være slået til (indstillingen anvender filtrene på din egen avatar og er slået til som standard), genindlæs avataren, og betragt den i et spejl.

## Relaterede sider [#related]

[Skalering og frasortering](/avatars/scaling-and-culling) beskriver, hvad der sker med dynamikken på andre spilleres avatarer, når de frasorteres. [CVR Avatar](/cck/components/cvr-avatar) er rodkomponenten, og [CVR Pointer](/cck/components/cvr-pointer) forklarer, hvorfor pointere ikke bør sidde under Magica Cloth.
