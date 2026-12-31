---
title: "Dynamik med Dynamic Bones, Magica Cloth och vind"
description: "Dynamic Bones, Magica Cloth 1 och 2 och vindzoner på avatarer och props i ChilloutVR: inbördes kollisioner, nätsynkad gravitation, teleportering, filter."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "e823aa84bea6"
---

Sekundär rörelse är allt som svänger, studsar eller fladdrar av sig självt, exempelvis hår, svansar, öron, kjolar och tyg. ChilloutVR använder tre system för detta, Dynamic Bones, Magica Cloth 1 och Magica Cloth 2. Här beskrivs hur spelet hanterar systemen när en avatar eller prop har lästs in, vilka inställningar för synlighetsgallring som åsidosätts, hur andra spelares händer påverkar dynamiken, hur vind och gravitation tillämpas och vad betraktarens innehållsfilter tar bort.

## System som stöds [#supported-systems]

Inget av de tre systemen ingår i CCK. Importera respektive paket från Unity Asset Store till projektet och använd komponenterna som vanligt. CCK har ingen tilläggsmodul för dem. Spelet har en egen kopia av varje system som används för att köra de sparade komponenterna.

| System | Tillåtet på | Anmärkning |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | avatarer, props, världar | Spelet använder en egen implementation, så vissa detaljer skiljer sig från versionen i Asset Store. Komponenter med flera rötter tillämpar fördelningskurvorna på varje rot. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | avatarer, props, världar | Mesh cloth, bone cloth och bone spring fungerar. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` och tillhörande colliders) | avatarer, props, världar | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` och vindkomponenterna i Magica Cloth 1 tillåts bara i världar. |
| Unitys `Cloth` | bara världar | Tas bort från avatarer och props. |

Magica Cloth 2 är en betald resurs som köps separat. Spelet refererar till den via det vanliga assemblynamnet `MagicaClothV2`, så importera paketet i originalskick och byt inte namn på assemblydefinitionen. Kontrollera i versionsanteckningarna vilken version av Magica Cloth 2 som ingår i spelet innan paketet i projektet uppdateras.

## Spelets inställningar för synlighetsgallring [#culling-settings-the-game-enforces]

När en avatar eller prop läses in skriver spelet över Magica-komponenternas inställningar för synlighetsgallring utifrån kameran. Värdena i Inspector gäller därför inte alltid i spelet.

| Komponent | Den egna avataren | Övriga kopior (andra spelares avatarer och alla props) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, mesh cloth | Camera Culling `Off` | Camera Culling `Keep` (paus medan tyget är dolt), metoden `ManualRenderer` med tygets egna källrenderare som underlag för synlighetsgallringen |
| Magica Cloth 2, bone cloth och bone spring | Camera Culling `Off` | De valda inställningarna behålls |
| Magica Cloth 1, alla typer av tyg | Synlighetsläget åsidosätts | Synlighetsläget åsidosätts för mesh cloth. För övriga typer behålls de valda inställningarna |

Tyget på den egna avataren pausas aldrig, så simuleringen fortsätter när spelaren tittar bort eller använder en spegel. Med standardläget `AnimatorLinkage` följer bone cloth i Magica Cloth 2 avatarens `Animator`. Spelet ställer in varje avatars `Animator`, även på andra spelares kopior, på Always Animate. Magica tolkar det som synlighetsläget `Off`, vilket gör att bone cloth på andra spelares avatarer fortsätter att simuleras även när ingen av renderarna är synlig. Synlighetsgallring utifrån avstånd, synfält och rang inaktiverar fortfarande hela avataren, inklusive tyget (se [Skalning och synlighetsbegränsning](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)).

På avatarer stänger spelet också av Magicas egen teleporteringshantering (i Magica Cloth 2 sätts `teleportMode` till läget för ingen hantering och i Magica Cloth 1 avmarkeras `ResetAfterTeleport`), eftersom spelet självt återställer tyget. Se [Teleportering](#teleports) nedan.

## Kollisioner mellan spelares innehåll [#intercollision]

Genom kollisioner mellan spelares innehåll kan en spelares colliders trycka undan en annan spelares Dynamic Bones och Magica Cloth 2. Varje betraktares inställningar under Settings > Interactions > Dynamic Bone Interaction styr detta helt, så funktionen kan inte tvingas på eller av från avataren. Magica Cloth 1 deltar inte.

| Inställning (nyckel) | Värden | Standardvärde | Funktion |
|---------------|--------|---------|------------------|
| Enable Interaction (`InteractionDynamicBoneInterCollisionEnabled`) | på, av | på | Huvudströmbrytare. |
| I can interact with (`InteractionDynamicBoneInterCollisionRelationFromMe`) | None, Friends, Everyone | Friends | Vilka spelares dynamik den lokala spelarens colliders får påverka. |
| Can interact with me (`InteractionDynamicBoneInterCollisionRelationForMe`) | None, Friends, Everyone | Friends | Vilka spelares colliders som får påverka den lokala spelarens dynamik. |
| Global Interaction (`InteractionDynamicBoneInterCollisionRelationGlobal`) | None, Friends, Everyone | None | Kollisioner mellan två andra parter. Med Friends måste båda vara vänner med den lokala spelaren. |
| Collision Placement (`InteractionDynamicBoneInterCollisionPlacement`) | Hands, HandAndFingers, Everything | Hands | Vilka colliders som delas, beroende på vilket humanoidben de sitter under. |

En colliders placering bestäms av det närmaste humanoidbenet uppåt i föräldrahierarkin (högst 20 nivåer bort). Hands delar colliders under höger eller vänster handben, HandAndFingers räknar också med fingerbenen och Everything delar alla colliders, även de som inte sitter under något humanoidben.

Spelet räknar bara avatarer som den lokala spelarens egna eller som vänners. Props får sin vänstatus från spelaren som spawnade dem. En prop som den lokala spelaren själv har spawnat räknas varken som egen eller som en väns. Med standardinställningen Friends påverkar den lokala spelarens händer därför inte tyget på spelarens egna props. För det krävs Everyone.

### Handcolliders som standard [#default-hand-colliders]

För att händerna ska fungera på alla humanoida avatarer lägger spelet till en Dynamic Bone-collider och en kapselcollider för Magica Cloth 2 på båda handbenen om ingen collider av respektive typ finns under handen. Storleken bestäms utifrån handbenens uppmätta längder. Om det redan finns en collider av rätt typ någonstans under handen används den och märks som handcollider i stället för att en ny läggs till. Egna handcolliders gör det möjligt att styra hur stora händerna upplevs när de påverkar andra spelares dynamik.

### Colliders som delas [#which-colliders-are-shared]

För Dynamic Bones undantas en collider om `Bound` är `Inside`, om den är en plancollider eller om storleken överstiger `0.5`. Storleken beräknas som den största skalningsfaktorn i världskoordinater multiplicerad med det största värdet av radien, den andra radien och höjden. För Magica Cloth 2 delas aldrig plancolliders.

En Dynamic Bone-collider kan hållas privat genom att ange `NIC` inom hakparenteser i dess GameObject-namn, exempelvis `HandCollider [NIC]`. När collidern startar gör spelet en skiftlägeskänslig matchning mot mönstret `\[.*NIC.*\]` och stänger av kollisioner mellan spelares innehåll för den. Collidern påverkar då fortfarande de egna benen, men inga andras. Det finns ingen motsvarande namnmärkning för Magica Cloth 2-colliders.

### Globala kollisioner i Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Sedan 2026.4.0 använder Magica Cloth 2 en gemensam pool av colliders för kollisioner mellan spelares innehåll, i stället för att lägga till varje tillåten collider på varje tyg. Varje tyg får bara colliders från avatarer och props vars referenspunkt ligger inom 3 m från tygets egen referenspunkt. Spelet uppdaterar poolen ungefär en gång i sekunden. Det förhindrar korta frysningar i välbesökta instanser där Global Interaction är aktiverat. Kollisioner mellan spelares Dynamic Bones har ingen sådan avståndsgräns.

## Vind [#wind]

En enda vindkälla i en prop eller värld räcker för alla system. Använd Unitys `WindZone` eller Magica Cloth 2-komponenten `MagicaWindZone` (vindkomponenterna i Magica Cloth 1 fungerar bara i världar). Vinden påverkar Unitys egen vind (terrängträd och allt annat som läser Unitys Wind Zones), Magica Cloth 1, Magica Cloth 2 och Dynamic Bones. När innehållet läses in lägger spelet till motsvarande vind för övriga system på samma objekt, med inställningarna i tabellen nedan. Vind från en Magica-komponent får dessutom Unitys vind att följa objektets rotation.

Vindkällor tillåts bara på props och i världar. Unity Wind Zones och `MagicaWindZone` är inte tillåtna på avatarer, så en avatar kan inte blåsa på sitt eget hår. Den tidigare vindinställningen för Dynamic Bones har tagits bort. Vind påverkar alltid Dynamic Bones, och betraktare kan ta bort vindzoner från props med innehållsfiltret Wind Zones.

| Placerad komponent | Resultat | Värden som kopieras från komponenten | Värden som inte kopieras |
|-----------|---------|----------------------------|------------|
| Unitys `WindZone`, Directional | Global directional | Main, Turbulence, Pulse Magnitude, Pulse Frequency. Riktningen följer objektets framåtriktning. | |
| Unitys `WindZone`, Spherical | Sphere radial | Main, Turbulence, Pulse Magnitude, Pulse Frequency | Radius. Zonen får alltid radien `10`, och spelet sätter även Unity-zonens Radius till `10`. |
| `MagicaWindZone` | Samma läge: global, sphere, box eller sphere radial | Main, turbulens, riktningsvinklar, dämpning, flaggan för additiv vind samt radie eller boxstorlek | Pulsstyrka och pulsfrekvens |
| Riktad vind i Magica Cloth 1 | Global directional | Main, turbulens, frekvens, riktning | Pulsstyrka |
| Områdesvind i Magica Cloth 1 | Box directional eller sphere directional | Main, turbulens, frekvens, riktning, områdets radie och storlek | Dämpning |

Värden som inte kopieras behåller spelets standardvärden. Styrkan är `5` (intervall `0` till `30`), turbulensen `1`, radien `10`, boxstorleken `10` längs varje axel, riktningsvinklarna `0`, pulsstyrkan `0.5` och pulsfrekvensen `0.5`. Dämpningskurvan avtar mjukt från `1` i mitten till `0` vid kanten, och vinden är inte additiv. Dynamic Bones beräknar radien för en sfärisk zon som zonens radie multiplicerad med objektets X-skala och mäter en boxzon i objektets lokala koordinater. Om objektet skalas ändras därför zonens storlek.

| Läge | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| Global directional | Directional | Global | Directional wind |
| Sphere directional | Directional | Sphere | Area wind med radien |
| Box directional | Directional | Box | Area wind med boxstorleken |
| Sphere radial | Spherical | Sphere radial | Area wind med radien |

### Kombination av vindzoner i Dynamic Bones [#how-dynamic-bones-combine-zones]

Dynamic Bones summerar vind på samma sätt som Magica Cloth 2. Varje bildruta samplar spelet vinden i en punkt per uppsättning Dynamic Bones (mittpunkten för avatarens eller propens ben), inte vid varje ben.

1. Räkna med varje zon som ger en märkbar kraft i punkten. En global zon räknas som oändligt stor.
2. Använd den zon med minst volym bland de icke-additiva zonerna som grundkraft. En liten zon med vindbyar i en världsomspännande vind ersätter därmed den större zonens vind.
3. Lägg till kraften från högst tre additiva zoner i den ordning de aktiverades. Ytterligare additiva zoner ignoreras.

## Gravitation [#gravity]

Gravitationszoner och ändrad gravitation i världen påverkar även dynamiken. Riktningen synkroniseras över nätverket. Spelarens klient skickar den gravitation som tillämpas på spelaren i rörelsedata, och alla andra klienter tillämpar riktningen på Dynamic Bones, Magica Cloth 1 och Magica Cloth 2 på sin kopia av avataren. Alla ser därför håret falla åt samma håll. Se [Gravity Zone](/cck/components/gravity-zone) för information om själva zonerna.

## Teleportering [#teleports]

Vid teleportering utan interpolering, exempelvis när spelaren spawnas igen, återställer både bärarens klient och alla andra klienter avatarens Dynamic Bones, Magica Cloth 1 och Magica Cloth 2 med bibehållen pose. Hår och tyg flyttas direkt till den nya positionen i stället för att sträckas ut över världen eller börja darra. Det är därför spelet stänger av Magicas egen teleporteringsdetektering på avatarer.

## Inaktivering av Dynamic Bones [#disabling-dynamic-bones]

När en `DynamicBone` som spelet redan simulerar inaktiveras, exempelvis av en animation som växlar komponenten eller dess GameObject, återställer spelet benens lokala positioner och rotationer till värdena från när komponenten konfigurerades. Rotbenet behåller sin position och får bara tillbaka sin rotation om det inte förgrenar sig i flera barn. Före build 27541677 (2026-12-20) behöll benen sin senaste simulerade pose.

## Innehållsfilter [#content-filters]

Betraktarens innehållsfilter kan ta bort dynamik från en avatar eller prop innan den visas. Varje post under Removables i Settings > Content Filters kan ställas in på Hide, Friends eller Show. Standardvärdena finns i [Innehållsfiltrering](/cck/content-filtering). Tabellen visar vad varje filter tar bort från dynamiksystemen.

| Filter | Tar bort |
|--------|---------|
| Bone Dynamics | `DynamicBone`, bone cloth och bone spring från Magica Cloth 2 samt `MagicaBoneCloth` och `MagicaBoneSpring` från Magica Cloth 1 |
| Cloth Dynamics | Mesh cloth från Magica Cloth 2 samt `MagicaMeshCloth` från Magica Cloth 1 |
| Bone Dynamics och Cloth Dynamics tillsammans | `MagicaMeshSpring`, `MagicaRenderDeformer` och `MagicaVirtualDeformer` från Magica Cloth 1 |
| Dynamics Colliders | `DynamicBoneCollider`, `DynamicBonePlaneCollider` och alla colliders från Magica Cloth 1 och 2 |
| Wind Zones (bara props) | Unitys `WindZone` och `MagicaWindZone`, inklusive den vind som spelet lade till för dem |

Före 2026.4.0 tog filtret Cloth Dynamics bara bort mesh cloth från Magica Cloth 2 när även Bone Dynamics filtrerades bort. Nu tar varje filter bort sin tygtyp oberoende av det andra.

Bygg avataren så att den fortfarande ser riktig ut när dynamiken tas bort. En kjol som bara ser ut som en kjol medan tyget simuleras ser trasig ut för betraktare som filtrerar bort det. Testa genom att ställa in Bone Dynamics och Cloth Dynamics på Hide och låta Filter Own Avatar vara aktiverat (det tillämpar filtren på den egna avataren och är på som standard). Ladda sedan om avataren och kontrollera utseendet i en spegel.

## Vidare läsning [#related]

[Skalning och synlighetsbegränsning](/avatars/scaling-and-culling) beskriver vad som händer med dynamiken på andra spelares avatarer när de döljs. [CVR Avatar](/cck/components/cvr-avatar) är rotkomponenten och [CVR Pointer](/cck/components/cvr-pointer) förklarar varför pekare inte bör placeras under Magica Cloth.
