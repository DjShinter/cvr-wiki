---
title: "Dynamik med Dynamic Bones, Magica Cloth och vind"
description: "Sekundär rörelse på avatarer och props i den aktuella spelbuilden, med Dynamic Bones, Magica Cloth 1 och 2, kollisioner mellan spelares innehåll, vind via CVRWindZone, nätverkssynkroniserad gravitation, återställning vid teleportering och innehållsfiltrering."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "40a9c2c6f8bf"
---

Sekundär rörelse är rörelse som uppstår när till exempel hår, svansar, öron, kjolar och tyg svänger, studsar eller fladdrar. ChilloutVR använder Dynamic Bones, Magica Cloth 1 och Magica Cloth 2. När en avatar eller prop läses in kan spelet ändra inställningarna för synlighetsbegränsning, koppla in kollisioner från andra spelares händer, tillämpa vind och gravitation och ta bort komponenter enligt betraktarens innehållsfilter.

## System som stöds [#supported-systems]

Inget av systemen ingår i CCK. Paketen importeras från Unity Asset Store och komponenterna används som vanligt, utan tilläggsmodul för CCK. Spelet använder en egen kopia av varje system för att köra de serialiserade komponenterna.

| System | Tillåtet på | Anmärkning |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | avatarer, props, världar | Spelet kör komponenterna i sin egen jobbaserade implementation (`Zettai.DbJobsAvatarManager`). Komponenter med flera rötter tillämpar fördelningskurvorna på varje rot. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | avatarer, props, världar | Stöds utan CCK-modul. Mesh cloth, bone cloth och bone spring fungerar. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` och tillhörande colliders) | avatarer, props, världar | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` och vindkomponenterna i Magica Cloth 1 tillåts bara i världar. |
| Unitys `Cloth` | bara världar | Tas bort från avatarer och props. |

Magica Cloth 2 köps separat. Spelet refererar till paketets vanliga assemblynamn `MagicaClothV2`, så paketet behöver importeras med sin ursprungliga assemblydefinition. Den aktuella spelbuilden anger inte vilken version av Magica Cloth 2 som ingår. Versionsanteckningarna anger vad som gäller inför en uppdatering av projektets kopia.

## Spelets inställningar för synlighetsbegränsning [#culling-settings-the-game-enforces]

När en avatar eller prop läses in ändrar spelet kamerans synlighetsinställningar på Magica-komponenterna. De värden som visas i Inspector gäller därför inte alltid i spelet.

| Komponent | Den egna avataren | Övriga kopior (andra spelares avatarer och alla props) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, mesh cloth | Camera Culling `Off` | Camera Culling `Keep` (paus medan tyget är dolt), metoden `ManualRenderer` och tygets egna källrenderare som underlag för synlighet |
| Magica Cloth 2, bone cloth och bone spring | Camera Culling `Off` | Inställningarna behålls |
| Magica Cloth 1, alla tyger | Synlighetsläget åsidosätts | Synlighetsläget åsidosätts för mesh cloth. Övriga inställningar behålls |

Tyget på den egna avataren fortsätter att simuleras när spelaren tittar bort eller använder en spegel. Med standardläget `AnimatorLinkage` följer bone cloth i Magica Cloth 2 avatarens `Animator`. Spelet ställer Animator på andra spelares avatarer till Cull Update Transforms, vilket motsvarar `Reset`. Därför återställs bone cloth när ingen av renderarna är synlig.

Spelet stänger också av Magicas egen teleporteringshantering på avatarer. I Magica Cloth 2 sätts `teleportMode` till läget för ingen hantering, och i Magica Cloth 1 stängs `ResetAfterTeleport` av. Spelet återställer tyget självt enligt avsnittet om [teleportering](#teleports).

## Kollisioner mellan spelares innehåll [#intercollision]

En spelares colliders kan påverka en annan spelares Dynamic Bones och Magica Cloth 2 genom kollisioner mellan spelares innehåll. `CVRDynamicsManager` hanterar kollisionerna helt enligt betraktarens inställningar, så de kan inte tvingas på eller av från avataren. Magica Cloth 1 deltar inte.

| Inställningsnyckel | Värden | Värde efter migrering av inställningar | Funktion |
|-------------|--------|-------------------------------------|------------------|
| `InteractionDynamicBoneInterCollisionEnabled` | på, av | på | Huvudströmbrytare. |
| `InteractionDynamicBoneInterCollisionRelationFromMe` | `None`, `Friends`, `Everyone` | `Friends` | Vilka spelares dynamik den lokala spelarens colliders får påverka. |
| `InteractionDynamicBoneInterCollisionRelationForMe` | `None`, `Friends`, `Everyone` | `Friends` | Vilka spelares colliders som får påverka den lokala spelarens dynamik. |
| `InteractionDynamicBoneInterCollisionRelationGlobal` | `None`, `Friends`, `Everyone` | `None` | Kollisioner mellan två andra parter. Med `Friends` måste båda vara vänner med den lokala spelaren. |
| `InteractionDynamicBoneInterCollisionPlacement` | `Hands`, `HandAndFingers`, `Everything` | `Hands` | Vilka colliders som delas, utifrån vilket humanoidben de sitter under. |

En colliders placering bestäms av närmaste humanoidben uppåt i hierarkin, högst 20 nivåer bort. `Hands` delar colliders under vänster eller höger handben. `HandAndFingers` räknar även med fingerbenen, medan `Everything` delar alla colliders, även de som inte sitter under något humanoidben.

Spelet betraktar bara spelares avatarer som den lokala spelarens egna eller som vänners. Props ärver vänstatus från spelaren som spawnade dem, men props som den lokala spelaren spawnade räknas varken som egna eller som vänners. Med standardvärdet `Friends` påverkar den lokala spelarens händer därför inte tyget på spelarens egna props. För det krävs `Everyone`.

### Förvalda handcolliders [#default-hand-colliders]

För att händerna ska fungera på alla humanoida avatarer lägger spelet till en Dynamic Bone-collider och en kapselcollider för Magica Cloth 2 på respektive handben om ingen collider av samma typ redan finns därunder. Storleken beräknas från handbenens längd. En befintlig collider av rätt typ under handen används och märks som handcollider. Egna handcolliders gör det därför möjligt att styra hur stor del av handen som påverkar andra spelares dynamik.

### Colliders som delas [#which-colliders-are-shared]

En collider för Dynamic Bones hoppas över om `Bound` är `Inside`, om den är plan eller om storleken överstiger `0.5`. Storleken beräknas genom att multiplicera den största skalningsfaktorn i världskoordinater med det största värdet av radien, den andra radien och höjden. Plana colliders för Magica Cloth 2 delas aldrig.

En Dynamic Bone-collider kan undantas från kollisioner med andra genom att skriva `NIC` inom hakparenteser i dess GameObject-namn, exempelvis `HandCollider [NIC]`. När collidern startar gör spelet en skiftlägeskänslig matchning mot `\[.*NIC.*\]` och stänger av delningen. Collidern påverkar fortfarande de egna benen. Magica Cloth 2 saknar motsvarande namnmärkning.

### Globala kollisioner i Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Sedan 2026.4.0 använder Magica Cloth 2 en gemensam pool för kollisioner mellan spelares innehåll. Tidigare lades alla tillåtna colliders till på varje tyg. Varje tyg får bara colliders från avatarer och props vars referenspunkt ligger inom 3 m från tygets referenspunkt. Poolen uppdateras ungefär en gång per sekund. Det minskar ryckigheten i välbesökta instanser där den globala relationen är aktiverad. Kollisioner mellan spelares Dynamic Bones har ingen sådan avståndsgräns.

## Vind [#wind]

All vind går genom `ABI.CCK.Components.CVRWindZone` i `Assembly-CSharp.dll`. Komponenten ingår inte i CCK. När en värld eller prop läses in lägger spelet till en `CVRWindZone` bredvid varje `WindZone` från Unity, `MagicaWindZone` från Magica Cloth 2 och vindkomponent från Magica Cloth 1. Spelet kopierar inställningarna dit och skapar motsvarande komponenter som saknas på samma objekt. En zon styr sedan både Unitys vind, till exempel för terrängträd och andra objekt som läser Unitys Wind Zone, och Magica Cloth 1 och 2 samt Dynamic Bones.

Vindkällor tillåts bara på props och i världar. Unitys Wind Zone, `MagicaWindZone` och `CVRWindZone` tas bort från avatarer, så en avatar kan inte blåsa på sitt eget hår. Den tidigare vindinställningen för Dynamic Bones har tagits bort och vind påverkar alltid Dynamic Bones. Vindzonsfiltret kan användas för att ta bort vindzoner från props.

| Fält i `CVRWindZone` | Standardvärde | Intervall | Anmärkning |
|---------------------|---------|-------|-------|
| `mode` | `GlobalDirectional` | | Se värdena nedan. |
| `windMain` | `5` | `0` till `30` | Styrka. |
| `windTurbulence` | `1` | `0` till `1` | |
| `radius` | `10` | | Sfäriska lägen. |
| `boxSize` | `(10, 10, 10)` | | Boxläge. |
| `directionAngleX`, `directionAngleY` | `0` | `-180` till `180` | Riktning relativt objektet för riktade lägen. |
| `windPulseMagnitude` | `0.5` | `0` till `1` | Skickas till Unitys vind. |
| `windPulseFrequency` | `0.5` | `0` till `10` | Skickas till Unitys vind och Magica Cloth 1. |
| `attenuation` | mjuk övergång från `1` till `0` | | Avtagande styrka från områdets mitt till kanten. |
| `isAddition` | `false` | | Additiv zon, se nedan. |

| Läge | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| `GlobalDirectional` | Directional | Global | `MagicaDirectionalWind` |
| `SphereDirectional` | Directional | Sphere | `MagicaAreaWind` med `radius` |
| `BoxDirectional` | Directional | Box | `MagicaAreaWind` med `boxSize` |
| `SphereRadial` | Spherical | Sphere radial | `MagicaAreaWind` med `radius` |

När befintliga komponenter konverteras blir Unitys Wind Zone i läget Directional till `GlobalDirectional`, medan läget Spherical blir `SphereRadial`. Styrkan, turbulensen och båda pulsvärdena behålls. En `MagicaWindZone` behåller läge, styrka, turbulens, riktning, dämpning, storlek och flaggan för additiv vind. Riktad vind i Magica Cloth 1 blir `GlobalDirectional` och områdesvind blir `BoxDirectional` eller `SphereDirectional`. Värden som saknas i källan får standardvärdena ovan.

### Kombination av vindzoner i Dynamic Bones [#how-dynamic-bones-combine-zones]

Dynamic Bones kombinerar vind på samma sätt som Magica Cloth 2. För varje bildruta läser spelet vinden i en punkt per uppsättning Dynamic Bones, vid mitten av avatarens eller propens ben.

1. Spelet räknar med varje zon som ger en märkbar kraft i punkten. En global zon räknas som oändligt stor.
2. Spelet använder den minsta icke-additiva zonen som grundkraft. En liten zon med vindbyar kan därför ersätta en kontinuerlig vind i hela världen.
3. Spelet lägger till kraften från högst tre additiva zoner i den ordning de aktiverades. Övriga additiva zoner ignoreras.

## Gravitation [#gravity]

Gravitationszoner och ändrad världsgravitation påverkar också dynamiken. Spelarens klient skickar den gravitationsriktning som tillämpas på spelaren i rörelsepaketet. Andra klienter tillämpar riktningen på Dynamic Bones, Magica Cloth 1 och Magica Cloth 2 på sina kopior av avataren. Klienterna behöver inte längre mäta gravitationen för varje avatar i instansen och alla ser håret falla åt samma håll. Se [Gravity Zone](/cck/components/gravity-zone) för information om zonerna.

## Teleportering [#teleports]

Vid teleportering utan interpolering, exempelvis vid respawn, ökar spelarens klient en kontinuitetsräknare i rörelsepaketet. Bärarens klient och alla andra klienter återställer då avatarens Dynamic Bones, Magica Cloth 1 och Magica Cloth 2 men behåller den aktuella posen. Hår och tyg flyttas direkt till den nya positionen utan att sträckas ut över världen eller börja darra. Därför stänger spelet av Magicas egen teleporteringsdetektering på avatarer.

## Innehållsfilter [#content-filters]

Betraktarens innehållsfilter kan ta bort dynamik innan en avatar eller prop visas. [Innehållsfiltrering](/cck/content-filtering) listar filtren och deras standardvärden. Tabellen visar vilka delar av dynamiksystemen de tar bort.

| Flagga i `Removable` | Tar bort |
|------------------|---------|
| `DynamicBones` | `DynamicBone`, bone cloth och bone spring från Magica Cloth 2 samt `MagicaBoneCloth` och `MagicaBoneSpring` från Magica Cloth 1 |
| `DynamicMesh` | Mesh cloth från Magica Cloth 2 samt `MagicaMeshCloth` från Magica Cloth 1 |
| `DynamicBones` och `DynamicMesh` tillsammans | `MagicaMeshSpring`, `MagicaRenderDeformer` och `MagicaVirtualDeformer` från Magica Cloth 1 |
| `DynamicsColliders` | `DynamicBoneCollider`, `DynamicBonePlaneCollider` och samtliga colliders från Magica Cloth 1 och 2 |
| `WindZone` | `WindZone` från Unity, `MagicaWindZone` och `CVRWindZone` på props |

Före 2026.4.0 tog filtret Dynamic Mesh bara bort mesh cloth från Magica Cloth 2 om även Dynamic Bones filtrerades bort. Nu tar varje filter bort sin tygtyp oberoende av det andra.

Avataren behöver se riktig ut även när dynamiken tas bort. En kjol som bara får sin form när tyget simuleras ser fel ut för betraktare som filtrerar bort det.

## Vidare läsning [#related]

[Skalning och synlighetsbegränsning](/avatars/scaling-and-culling) beskriver vad som händer med dynamiken när andra spelares avatarer döljs. [CVR Avatar](/cck/components/cvr-avatar) är rotkomponenten och [CVR Pointer](/cck/components/cvr-pointer) beskriver varför pekare bör placeras utanför Magica Cloths hierarki.
